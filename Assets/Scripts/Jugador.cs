using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    /// <summary>
    /// Bici arcade: pedalea, gira, se pega a rampas y cuartos de tubo, salta (con carga), hace giros,
    /// mortales y poses en el aire, grind en barandales, manual en el suelo y encadena combos.
    /// Aterrizar chueco, chocar de frente o contra un auto = caída.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Jugador : MonoBehaviour
    {
        public enum Estado { Normal, Grind, Caido, Estacionado }

        // ---------------------------------------------------------- estadísticas (las pone Juego según bici y accesorios)
        public float velMax = 12f, acel = 4.2f, saltoF = 1f, giroF = 1f, trucosF = 1f, tolerancia = 38f, agarre = 1f, amortiguacion;
        public float turbo; // segundos restantes de turbo
        float enRampa;                 // >0: acabamos de subir una rampa con el potenciador
        public float ImpulsoVisual;    // para el destello "IMPULSO" del HUD
        public float Equilibrio;       // -1..1 en un agarre de barra (0 = centrado)
        public bool EnAgarre => estado == Estado.Grind;

        // ---------------------------------------------------------- estado público
        public Estado estado = Estado.Normal;
        public bool EnSuelo { get; private set; }
        public float Velocidad => velocidad;
        public Vector3 Adelante => adelante;
        public Vector3 AdelantePlano { get { var a = adelante; a.y = 0; return a.sqrMagnitude > .001f ? a.normalized : transform.forward; } }
        public float TiempoAire => tiempoAire;
        public int ComboPuntos => comboPuntos;
        public int ComboMult => comboMult;
        public string ComboTexto => comboTexto;
        public float CargaSalto => carga;
        public bool EnManual => enManual;
        public float DistanciaRecorrida;

        Rigidbody rb;
        float velocidad, tiempoAire, tiempoDesdeSalto = 1f, carga;
        Vector3 adelante = Vector3.forward, normal = Vector3.up, despegueNormal = Vector3.up;
        bool vertAire;
        float giroAcum, mortalAcum, poseTiempo, giroVisualVert;
        float giroObj, mortalObj, barspin, barspinObj, poseT, manualT;
        string poseNombre = "Superman";
        bool poseActiva, poseUsada;
        float fuerzaSalto;
        bool biciMeshy;
        Brecha brechaPendiente;
        float velAnterior;

        // combo
        int comboPuntos, comboMult;
        string comboTexto = "";
        float comboTimer;
        bool comboVivo;
        readonly List<string> trucosCombo = new List<string>();

        // grind
        Riel riel;
        float sRiel, dirRiel, enfriarRiel;
        Riel rielAnterior;
        float tiempoGrind;

        // manual
        bool enManual;
        float tiempoManual;

        // caída
        float timerCaida;

        // visual
        public Transform pivote;
        public BiciVisual bici;
        public CiclistaVisual ciclista;
        public Jinete jinete;
        Light faro;
        float anguloRuedas, anguloBielas, inclinacion, direccionVisual;
        float bamboleo;

        const float AlturaPivote = .75f;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.mass = 80f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.freezeRotation = true;
            rb.useGravity = true;
            rb.linearDamping = 0f;
            gameObject.layer = 2; // Ignore Raycast: los rayos de la bici no se ven a sí mismos
            var s1 = gameObject.AddComponent<SphereCollider>();
            s1.center = new Vector3(0, .75f, -.1f); s1.radius = .42f;
            var s2 = gameObject.AddComponent<SphereCollider>();
            s2.center = new Vector3(0, .75f, .55f); s2.radius = .25f;
            var mat = new PhysicsMaterial("Bici") { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum, bounciness = 0f };
            s1.sharedMaterial = mat; s2.sharedMaterial = mat;

            pivote = new GameObject("Pivote").transform;
            pivote.SetParent(transform, false);
            pivote.localPosition = new Vector3(0, AlturaPivote, 0);

            var luz = new GameObject("FaroLuz");
            faro = luz.AddComponent<Light>();
            faro.type = LightType.Spot;
            faro.spotAngle = 55f;
            faro.range = 18f;
            faro.intensity = 2.2f;
            faro.color = new Color(1f, .96f, .88f);
            faro.shadows = LightShadows.None;
            faro.renderMode = LightRenderMode.ForcePixel;
            faro.enabled = false;
        }

        // ---------------------------------------------------------- apariencia

        public void Vestir(Articulo tipoBici, Color colorBici, Atuendo atuendo)
        {
            for (int i = pivote.childCount - 1; i >= 0; i--) Destroy(pivote.GetChild(i).gameObject);
            var cont = new GameObject("Modelo").transform;
            cont.SetParent(pivote, false);
            cont.localPosition = new Vector3(0, -AlturaPivote, 0);
            bici = Modelos.Bici(tipoBici, colorBici, cont);
            ciclista = Modelos.Ciclista(atuendo, bici, cont);
            // bici de Meshy si existe: se ocultan las piezas hechas por código (las piernas siguen pedaleando)
            string f = tipoBici != null ? tipoBici.forma : "urbana";
            string meshy = f == "bmx" ? "bici-bmx" : (f == "montana" || f == "fat" ? "bici-montana" : (f == "carreras" ? "bici-ruta" : "bici-urbana"));
            biciMeshy = ModelosForja.Tiene(meshy);
            if (biciMeshy)
            {
                foreach (var r in bici.raiz.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                float largo = f == "bmx" ? 1.55f : (f == "fat" ? 1.85f : 1.75f);
                var go = ModelosForja.Objeto(meshy, bici.raiz, largo, false, colorBici, true, false, true);
                if (go != null && f == "fat") go.transform.localScale = new Vector3(1.4f, 1f, 1f);
            }
            // repartidor de Meshy montado (IK a pedales y manubrio); si no existe, queda el hecho por código
            jinete = Jinete.Crear(ciclista.raiz, bici, atuendo);
            if (jinete != null)
                foreach (var r in ciclista.raiz.GetComponentsInChildren<Renderer>(true))
                    if (!r.transform.IsChildOf(jinete.modelo)) r.enabled = false;
            Sombras.Agregar(cont.gameObject);
            faro.transform.SetParent(bici.faro, false);
            faro.transform.localPosition = Vector3.zero;
            faro.transform.localRotation = Quaternion.Euler(8, 0, 0);
        }

        /// <summary>Bici estacionada para las escenas a pie: quieta y sin ciclista.</summary>
        public void Estacionar(bool si)
        {
            if (si)
            {
                if (estado == Estado.Grind || estado == Estado.Caido) Levantarse();
                estado = Estado.Estacionado;
                rb.linearVelocity = Vector3.zero;
                rb.isKinematic = true;
                velocidad = 0;
                PerderCombo(false);
                ReiniciarAire();
                pivote.localRotation = Quaternion.Euler(0, 0, 9f); // apoyada en la pata
            }
            else
            {
                rb.isKinematic = false;
                estado = Estado.Normal;
                pivote.localRotation = Quaternion.identity;
            }
            if (ciclista != null) ciclista.raiz.gameObject.SetActive(!si);
        }

        public void ConfigurarFaro(bool noche, float alcance)
        {
            faro.enabled = noche;
            faro.range = alcance;
            faro.intensity = alcance > 40 ? 3f : 2.2f;
        }

        public void Reaparecer(Vector3 pos, Vector3 dir)
        {
            estado = Estado.Normal;
            transform.position = pos + Vector3.up * .3f;
            rb.position = transform.position;
            rb.linearVelocity = Vector3.zero;
            dir.y = 0;
            adelante = dir.sqrMagnitude > .01f ? dir.normalized : Vector3.forward;
            normal = Vector3.up;
            velocidad = 0;
            EnSuelo = false;
            ReiniciarAire();
            PerderCombo(false);
            pivote.localRotation = Quaternion.identity;
            if (ciclista != null) ciclista.raiz.localPosition = Vector3.zero;
            rb.rotation = Quaternion.LookRotation(adelante);
        }

        public void Frenar(float factor) { velocidad *= factor; rb.linearVelocity *= factor; }

        // ---------------------------------------------------------- física

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            fuerzaSalto = Controles.SaltoFuerza;
            Controles.SaltoFuerza = 0;
            bool soltoSalto = fuerzaSalto > 0;
            if (estado == Estado.Estacionado) return;
            if (turbo > 0) turbo -= dt;
            if (enRampa > 0) enRampa -= dt;
            if (ImpulsoVisual > 0) ImpulsoVisual -= dt * 1.5f;
            if (enfriarRiel > 0) enfriarRiel -= dt;

            if (estado == Estado.Caido)
            {
                timerCaida -= dt;
                rb.linearVelocity = new Vector3(rb.linearVelocity.x * .92f, rb.linearVelocity.y, rb.linearVelocity.z * .92f);
                if (timerCaida <= 0) Levantarse();
                return;
            }
            if (estado == Estado.Grind) { PasoGrind(dt, soltoSalto); velAnterior = velocidad; return; }

            tiempoDesdeSalto += dt;
            Vector3 arriba = EnSuelo ? normal : Vector3.up;
            Vector3 origen = rb.position + arriba * .9f;
            bool toca = Physics.SphereCast(origen, .22f, -arriba, out RaycastHit h, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float altura = toca ? h.distance + .22f - .9f : 99f;
            bool suelo = toca && tiempoDesdeSalto > .15f && h.normal.y > -.3f &&
                         (EnSuelo ? altura < .55f : (altura < .18f && Vector3.Dot(rb.linearVelocity, h.normal) < 1.5f));
            if (EnSuelo && toca && Vector3.Angle(h.normal, normal) > 50f && altura > .1f) suelo = false; // borde brusco: despega

            if (suelo)
            {
                if (!EnSuelo) Aterrizar(h.normal);
                if (estado == Estado.Caido) return;
                EnSuelo = true;
                normal = Vector3.Slerp(normal, h.normal, .6f).normalized;
                PasoSuelo(dt, altura, soltoSalto);
            }
            else
            {
                if (EnSuelo) Despegar();
                EnSuelo = false;
                PasoAire(dt);
            }
            velAnterior = velocidad;
            DistanciaRecorrida += rb.linearVelocity.magnitude * dt;
        }

        float VelObjetivo()
        {
            float f = Juego.Instancia != null ? Juego.Instancia.FactorAgua : 1f;
            float s = Juego.Instancia != null ? Juego.Instancia.FactorSalud : 1f;
            return velMax * f * s * (turbo > 0 ? 1.3f : 1f);
        }

        void PasoSuelo(float dt, float altura, bool soltoSalto)
        {
            // velocidad real (los choques la reducen)
            Vector3 proy = Vector3.ProjectOnPlane(adelante, normal);
            if (proy.sqrMagnitude > .0004f) adelante = proy.normalized;
            velocidad = Vector3.Dot(rb.linearVelocity, adelante);

            float objetivo = VelObjetivo();
            // pedales: el ritmo (alternar izquierdo y derecho) fija la velocidad meta
            float pedal = Controles.Pedal * (Juego.Instancia != null ? Juego.Instancia.FactorEnergia : 1f);
            if (Controles.Freno) velocidad = Mathf.MoveTowards(velocidad, 0f, 10f * Clima.Agarre * dt);
            else if (pedal > .02f)
            {
                float meta = objetivo * Mathf.Clamp01(.2f + pedal * .9f);
                if (velocidad < meta) velocidad += acel * (.4f + pedal) * Mathf.Sqrt(Mathf.Clamp01(1f - velocidad / Mathf.Max(.1f, meta)) + .05f) * dt;
                else velocidad = Mathf.MoveTowards(velocidad, meta, .8f * dt);
            }
            velocidad -= velocidad * .06f * dt;
            // pendientes. En rampas: potenciador que no deja que la gravedad te regrese y te lleva a la
            // velocidad de salto (más alta mientras más empinada); al despegar suma un impulso hacia arriba
            float subida = -Vector3.Dot(Physics.gravity, adelante);
            if (subida > 1.2f && velocidad > .8f && !Controles.Freno && normal.y < .985f)
            {
                float minimo = Mathf.Lerp(9f, 13.5f, Mathf.InverseLerp(1.2f, 7f, subida));
                if (velocidad < minimo) velocidad = Mathf.MoveTowards(velocidad, minimo, 22f * dt);
                enRampa = .3f;
                ImpulsoVisual = 1f;
                if (turbo < .5f) turbo = .5f;
            }
            else velocidad += Vector3.Dot(Physics.gravity, adelante) * dt * .9f;
            velocidad = Mathf.Clamp(velocidad, -3f, 34f);

            // girar alrededor de la normal
            float v = Mathf.Abs(velocidad);
            float tasa = Mathf.Lerp(150f, 70f, v / 16f) * giroF * agarre * Clima.Agarre;
            if (v < .5f) tasa = 95f;
            adelante = Quaternion.AngleAxis(Controles.Giro * tasa * dt, normal) * adelante;

            // manual (caballito): mantiene vivo el combo
            while (Controles.SacarGesto(out Gesto gs))
                if (gs == Gesto.Arriba || gs == Gesto.Abajo) manualT = 2.6f;
            if (manualT > 0) manualT -= dt;
            if (manualT > 0 && velocidad > 2.5f && normal.y > .8f)
            {
                if (!enManual) { enManual = true; tiempoManual = 0; AgregarTruco("Manual", 150); }
                tiempoManual += dt;
                comboPuntos += Mathf.RoundToInt(80 * dt * 10) / 10;
                comboTimer = 1.3f;
            }
            else enManual = false;

            // salto (movimiento brusco del teléfono hacia arriba)
            if (soltoSalto)
            {
                carga = fuerzaSalto;
                float imp = (4.3f + 3.2f * fuerzaSalto) * saltoF;
                rb.linearVelocity = adelante * velocidad + normal * imp;
                carga = 0;
                EnSuelo = false;
                tiempoDesdeSalto = 0;
                Despegar();
                Sonidos.Reproducir("salto", .5f);
                return;
            }

            // pegarse a la superficie
            float corr = Mathf.Clamp(-altura * 12f, -6f, 3f);
            rb.linearVelocity = adelante * velocidad + normal * (corr - .5f);
            rb.MoveRotation(Quaternion.LookRotation(adelante, normal));

            // combo: se cierra si pasa tiempo en el suelo sin trucos
            if (comboVivo && !enManual)
            {
                comboTimer -= dt;
                if (comboTimer <= 0) CerrarCombo();
            }
        }

        void Despegar()
        {
            tiempoAire = 0;
            despegueNormal = normal;
            vertAire = normal.y < .45f && Vector3.Dot(rb.linearVelocity, Vector3.up) > 1f;
            if (vertAire)
            {
                // salida de cuarto de tubo: sube recto y regresa a la rampa
                Vector3 plano = new Vector3(normal.x, 0, normal.z).normalized;
                float sube = Mathf.Max(rb.linearVelocity.magnitude, 3f);
                rb.linearVelocity = Vector3.up * sube + plano * .35f;
                giroVisualVert = 0;
            }
            else if (enRampa > 0)
            {
                // salida de rampa con potenciador: salto alto y largo en cualquier rampa
                rb.linearVelocity += (normal * 2.4f + Vector3.up * 1.8f) * saltoF;
                enRampa = 0;
                Sonidos.Reproducir("salto", .6f);
            }
            enManual = false;
        }

        void PasoAire(float dt)
        {
            tiempoAire += dt;
            rb.AddForce(Physics.gravity * .45f, ForceMode.Acceleration);

            Vector3 plano = new Vector3(adelante.x, 0, adelante.z);
            if (plano.sqrMagnitude < .01f) plano = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
            if (plano.sqrMagnitude < .01f) plano = transform.forward;
            plano.Normalize();
            if (!vertAire) plano = Quaternion.AngleAxis(Controles.Giro * 70f * dt, Vector3.up) * plano;
            adelante = Vector3.Slerp(adelante, plano, 4f * dt).normalized;
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, Quaternion.LookRotation(plano, Vector3.up), 5f * dt));

            if (vertAire) giroVisualVert = Mathf.MoveTowards(giroVisualVert, 180f, 260f * dt);

            // trucos
            // trucos con gestos: cada gesto pide una vuelta completa que se va haciendo en el aire
            while (Controles.SacarGesto(out Gesto g))
            {
                switch (g)
                {
                    case Gesto.Arriba: mortalObj += 360f; break;
                    case Gesto.Abajo: mortalObj -= 360f; break;
                    case Gesto.Derecha: giroObj += 360f; break;
                    case Gesto.Izquierda: giroObj -= 360f; break;
                    case Gesto.DosDedos: barspinObj += 360f; break;
                    case Gesto.Pellizcar: poseNombre = "Sin manos"; poseT = .8f; break;
                    case Gesto.Abrir: poseNombre = "Superman"; poseT = .95f; break;
                }
            }
            giroAcum = Mathf.MoveTowards(giroAcum, giroObj, 640f * trucosF * dt);
            mortalAcum = Mathf.MoveTowards(mortalAcum, mortalObj, 470f * trucosF * dt);
            barspin = Mathf.MoveTowards(barspin, barspinObj, 1000f * trucosF * dt);
            if (poseT > 0) { poseT -= dt; poseActiva = true; poseUsada = true; poseTiempo += dt; }
            else if (Controles.Manteniendo) { poseNombre = "Can-can"; poseActiva = true; poseUsada = true; poseTiempo += dt; }
            else poseActiva = false;
            carga = 0;

            // brechas
            if (brechaPendiente == null)
            {
                Vector3 c = rb.position + Vector3.up * .8f;
                foreach (var b in Mundo.brechas) if (b.Contiene(c)) { brechaPendiente = b; break; }
            }

            // grind al caer sobre un barandal
            if (rb.linearVelocity.y < 1.5f && Mundo.rieles.Count > 0) BuscarRiel();
        }

        void BuscarRiel()
        {
            Vector3 p = rb.position;
            Vector3 vh = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
            if (vh.magnitude < 2f) return;
            foreach (var r in Mundo.rieles)
            {
                if (r == rielAnterior && enfriarRiel > 0) continue;
                Vector3 q = Geometria.CercanoSegmento(p, r.a, r.b, out float t);
                Vector3 d = p - q;
                // si saltaste hace poco, la bici "se agarra" de barras más altas o algo alejadas
                bool salto = tiempoDesdeSalto < 1.8f;
                float tolY = salto ? 1.35f : .55f, tolH = salto ? 1.1f : .6f;
                if (d.y > .55f || d.y < -tolY || new Vector2(d.x, d.z).magnitude > tolH) continue;
                Vector3 dirR = r.Dir;
                float alineado = Vector3.Dot(vh.normalized, new Vector3(dirR.x, 0, dirR.z).normalized);
                if (Mathf.Abs(alineado) < (salto ? .4f : .55f)) continue;
                if ((t <= .01f && alineado < 0) || (t >= .99f && alineado > 0)) continue;
                EmpezarGrind(r, t, alineado > 0 ? 1f : -1f, vh.magnitude);
                return;
            }
        }

        void EmpezarGrind(Riel r, float t, float dir, float rapidez)
        {
            // un grind también es aterrizar: valida los trucos del aire
            if (!ValidarTrucosAire(true)) return;
            estado = Estado.Grind;
            riel = r; sRiel = t * r.Largo; dirRiel = dir;
            velocidad = Mathf.Max(rapidez, 4f);
            tiempoGrind = 0;
            Equilibrio = Random.Range(-.18f, .18f);
            EnSuelo = false;
            AgregarTruco("Grind", 200);
            Sonidos.Reproducir("grind", .6f);
        }

        void PasoGrind(float dt, bool soltoSalto)
        {
            tiempoGrind += dt;
            velocidad = Mathf.Max(3f, velocidad - .8f * dt + Vector3.Dot(Physics.gravity, riel.Dir * dirRiel) * dt * .6f);
            sRiel += velocidad * dirRiel * dt;
            // barra de equilibrio: se inclina sola (cada vez más) y tú la corriges girando el teléfono
            float inestable = .9f + tiempoGrind * .1f;
            Equilibrio += (Equilibrio * inestable + (Mathf.PerlinNoise(Time.time * 1.4f, 7.3f) - .5f) * 1.7f) * dt;
            Equilibrio += Controles.Giro * 2.1f * dt;
            if (Mathf.Abs(Equilibrio) >= 1f)
            {
                estado = Estado.Normal;
                rielAnterior = riel; enfriarRiel = .6f;
                rb.linearVelocity = riel.Dir * dirRiel * velocidad * .5f + Vector3.up;
                riel = null;
                Equilibrio = 0;
                Caer("Perdiste el equilibrio en la barra");
                return;
            }
            float centrado = 1f - Mathf.Abs(Equilibrio);
            comboPuntos += Mathf.RoundToInt(120 * dt * 10 * (1f + centrado)) / 10 + 1;
            comboTimer = 1.3f;
            Vector3 dir = riel.Dir * dirRiel;
            Vector3 p = riel.a + riel.Dir * Mathf.Clamp(sRiel, 0, riel.Largo);
            rb.MovePosition(p + Vector3.up * .02f);
            rb.linearVelocity = dir * velocidad;
            adelante = dir;
            rb.MoveRotation(Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z).normalized, Vector3.up) * Quaternion.Euler(0, 0, -Equilibrio * 28f));
            bool fin = sRiel < 0 || sRiel > riel.Largo;
            if (fin || soltoSalto)
            {
                estado = Estado.Normal;
                rielAnterior = riel; enfriarRiel = .4f;
                Juego.Instancia?.RegistrarGrind(tiempoGrind * velocidad);
                rb.linearVelocity = dir * velocidad + Vector3.up * (soltoSalto ? 5f * saltoF : 1f);
                tiempoDesdeSalto = 0;
                riel = null;
                Despegar();
            }
        }

        /// <summary>Revisa los giros, mortales y poses al tocar suelo o riel. Devuelve false si te caes.</summary>
        bool ValidarTrucosAire(bool enRiel)
        {
            float tol = tolerancia;
            float devGiro = Mathf.Abs(Mathf.DeltaAngle(0, giroAcum));
            float devMortal = Mathf.Abs(Mathf.DeltaAngle(0, mortalAcum));
            string motivo = null;
            if (poseActiva) motivo = "¡Aterrizaste en pose!";
            else if (devGiro > tol * 1.3f) motivo = "¡Giro incompleto!";
            else if (devMortal > tol) motivo = "¡Mortal incompleto!";
            else if (Mathf.Abs(Mathf.DeltaAngle(0, barspin)) > 70f) motivo = "¡Barspin incompleto!";
            if (motivo != null) { Caer(motivo); return false; }

            int giros = Mathf.RoundToInt(Mathf.Abs(giroAcum) / 360f);
            int mortales = Mathf.RoundToInt(Mathf.Abs(mortalAcum) / 360f);
            int barspins = Mathf.RoundToInt(barspin / 360f);
            bool adelanteMortal = mortalAcum < 0;
            if (giros == 1) AgregarTruco("360", 500);
            else if (giros == 2) AgregarTruco("720", 1500);
            else if (giros >= 3) AgregarTruco(giros * 360 + "", 1000 * giros * giros / 3);
            if (mortales == 1) AgregarTruco(adelanteMortal ? "Mortal adelante" : "Mortal atrás", adelanteMortal ? 1300 : 1000);
            else if (mortales >= 2) AgregarTruco((mortales == 2 ? "Doble mortal" : "Triple mortal") + (adelanteMortal ? " adelante" : ""), 3000 * (mortales - 1));
            if (barspins > 0) AgregarTruco(barspins == 1 ? "Barspin" : "Barspin x" + barspins, 600 * barspins);
            if (poseUsada) AgregarTruco(poseNombre, 300 + Mathf.RoundToInt(poseTiempo * 400));
            if (tiempoAire > 1.1f && !enRiel) AgregarTruco("Aire grande", Mathf.RoundToInt(tiempoAire * 180));
            if (brechaPendiente != null)
            {
                AgregarTruco(brechaPendiente.nombre, brechaPendiente.puntos);
                Juego.Instancia?.BrechaSuperada(brechaPendiente, comboPuntos);
            }
            Juego.Instancia?.RegistrarAire(giros, mortales, poseUsada, tiempoAire);
            ReiniciarAire();
            return true;
        }

        void ReiniciarAire()
        {
            giroAcum = mortalAcum = poseTiempo = giroVisualVert = 0;
            giroObj = mortalObj = barspin = barspinObj = poseT = 0;
            poseActiva = poseUsada = false;
            brechaPendiente = null;
            vertAire = false;
            tiempoAire = 0;
        }

        void Aterrizar(Vector3 n)
        {
            bool grande = tiempoAire > .25f || Mathf.Abs(giroAcum) > 30 || Mathf.Abs(mortalAcum) > 30 || poseUsada || Mathf.Abs(barspin) > 30;
            float impacto = -Vector3.Dot(rb.linearVelocity, n);
            bool vert = vertAire;
            if (grande)
            {
                if (!ValidarTrucosAire(false)) return;
                float limite = 17f + amortiguacion * 12f;
                if (impacto > limite) { Caer("¡Caída demasiado alta!"); return; }
                if (impacto > 10f) Juego.Instancia?.DanarPaquete((impacto - 10f) * 2.2f * (1f - amortiguacion), false);
                Sonidos.Reproducir("aterrizar", Mathf.Clamp01(impacto / 14f));
            }
            else ReiniciarAire();

            if (vert)
            {
                Vector3 baja = Vector3.ProjectOnPlane(Vector3.down, n);
                adelante = baja.sqrMagnitude > .01f ? baja.normalized : -adelante;
            }
            else
            {
                Vector3 pr = Vector3.ProjectOnPlane(adelante, n);
                if (pr.sqrMagnitude > .001f) adelante = pr.normalized;
            }
            velocidad = Mathf.Max(0, Vector3.Dot(rb.linearVelocity, adelante)) * .97f;
            if (vert) velocidad = Mathf.Max(velocidad, rb.linearVelocity.magnitude * .9f);
            normal = n;
            comboTimer = 1.3f;
        }

        // ---------------------------------------------------------- combos

        void AgregarTruco(string nombre, int puntos)
        {
            comboVivo = true;
            comboPuntos += puntos;
            comboMult++;
            trucosCombo.Add(nombre);
            comboTexto = trucosCombo.Count > 4 ? "… + " + string.Join(" + ", trucosCombo.GetRange(trucosCombo.Count - 4, 4)) : string.Join(" + ", trucosCombo);
            comboTimer = 1.3f;
        }

        void CerrarCombo()
        {
            if (comboVivo && comboPuntos > 0)
            {
                int total = comboPuntos * Mathf.Max(1, comboMult);
                Juego.Instancia?.SumarPuntos(total, comboTexto, comboMult);
            }
            comboVivo = false; comboPuntos = 0; comboMult = 0; comboTexto = ""; trucosCombo.Clear();
        }

        void PerderCombo(bool avisar)
        {
            if (avisar && comboVivo && comboPuntos > 0) Juego.Instancia?.Notificar("Combo perdido", new Color(1f, .4f, .3f));
            comboVivo = false; comboPuntos = 0; comboMult = 0; comboTexto = ""; trucosCombo.Clear();
        }

        // ---------------------------------------------------------- caídas y choques

        public void Caer(string motivo)
        {
            if (estado == Estado.Caido) return;
            estado = Estado.Caido;
            timerCaida = 2.3f;
            PerderCombo(true);
            ReiniciarAire();
            riel = null;
            enManual = false;
            velocidad = 0;
            Juego.Instancia?.Caida(motivo, Mathf.Clamp(8f + velAnterior * 1.7f + (motivo.Contains("tren") ? 40f : 0f), 10f, 70f));
            Sonidos.Reproducir("choque", 1f);
        }

        void Levantarse()
        {
            estado = Estado.Normal;
            pivote.localRotation = Quaternion.identity;
            if (ciclista != null) { ciclista.raiz.localPosition = Vector3.zero; ciclista.raiz.localRotation = Quaternion.identity; }
            rb.linearVelocity = Vector3.zero;
            velocidad = 0;
            normal = Vector3.up;
            Vector3 p = rb.position;
            if (p.y < -2f || Physics.CheckSphere(p + Vector3.up * .8f, .3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                Juego.Instancia?.ReaparecerEnCalle();
        }

        void OnCollisionEnter(Collision c)
        {
            if (estado == Estado.Caido) return;
            if (c.collider.GetComponentInParent<Tren>() != null) { Caer("¡Te alcanzó el tren!"); return; }
            var auto = c.collider.GetComponentInParent<Vehiculo>();
            if (auto != null)
            {
                float rel = c.relativeVelocity.magnitude;
                if (rel > 6f || auto.Velocidad > 4f)
                {
                    auto.Golpeado(this);
                    Caer(auto.Persiguiendo ? "¡Te atraparon!" : "¡Choque con un auto!");
                }
                return;
            }
            if (c.contactCount == 0) return;
            Vector3 n = c.GetContact(0).normal;
            float frontal = -Vector3.Dot(n, AdelantePlano);
            if (frontal > .75f && Mathf.Abs(n.y) < .5f && velAnterior > 9.5f) Caer("¡Contra la pared!");
        }

        // ---------------------------------------------------------- visual

        void Update()
        {
            if (bici == null || estado == Estado.Estacionado) return;
            float dt = Time.deltaTime;
            if (estado == Estado.Caido)
            {
                pivote.localRotation = Quaternion.Slerp(pivote.localRotation, Quaternion.Euler(0, 0, 85), 8f * dt);
                if (ciclista != null)
                {
                    ciclista.raiz.localPosition = Vector3.Lerp(ciclista.raiz.localPosition, new Vector3(-.9f, -.3f, .6f), 5f * dt);
                    ciclista.raiz.localRotation = Quaternion.Slerp(ciclista.raiz.localRotation, Quaternion.Euler(10, 30, 70), 5f * dt);
                }
                return;
            }
            float v = estado == Estado.Grind ? velocidad : velocidad;
            anguloRuedas += v / Mathf.Max(.2f, bici.radio) * Mathf.Rad2Deg * dt;
            bici.ruedaDel.localRotation = Quaternion.Euler(anguloRuedas, 0, 0);
            bici.ruedaTras.localRotation = Quaternion.Euler(anguloRuedas, 0, 0);
            bool pedalea = EnSuelo && Controles.Pedal > 0 && velocidad < VelObjetivo() * .98f;
            anguloBielas += (pedalea ? Mathf.Max(220f, v * 32f) : (EnSuelo ? 0 : 60f)) * dt;
            bici.bielas.localRotation = Quaternion.Euler(anguloBielas, 0, 0);
            direccionVisual = Mathf.Lerp(direccionVisual, EnSuelo ? Controles.Giro * 22f : 0, 10f * dt);
            bici.manubrio.localRotation = Quaternion.Euler(0, direccionVisual, 0);

            // piernas a los pedales
            if (ciclista != null)
            {
                float a = anguloBielas * Mathf.Deg2Rad;
                Vector3 e = bici.eje;
                Vector3 pd = e + new Vector3(.14f, -Mathf.Cos(a) * .17f, Mathf.Sin(a) * .17f) + new Vector3(0, .04f, 0);
                Vector3 pi = e + new Vector3(-.14f, Mathf.Cos(a) * .17f, -Mathf.Sin(a) * .17f) + new Vector3(0, .04f, 0);
                Vector3 c = ciclista.cadera;
                if (enManual || (!EnSuelo && poseActiva)) c += new Vector3(0, .05f, -.15f);
                Modelos.Pierna(ciclista.musloD, ciclista.espinillaD, c + new Vector3(.1f, 0, 0), pd);
                Modelos.Pierna(ciclista.musloI, ciclista.espinillaI, c + new Vector3(-.1f, 0, 0), pi);
                if (jinete != null)
                {
                    bool sueltaPies = poseActiva && poseNombre != "Sin manos";
                    bool sueltaManos = poseActiva && poseNombre != "Can-can";
                    jinete.Actualizar(pi, pd, sueltaPies, sueltaManos, dt);
                }
            }

            // inclinación, trucos y manual
            float incl = EnSuelo ? -Controles.Giro * Mathf.Lerp(0, 24f, Mathf.Abs(velocidad) / 13f) : 0;
            inclinacion = Mathf.Lerp(inclinacion, incl, 6f * dt);
            bamboleo = Mathf.Lerp(bamboleo, enManual ? -24f + Mathf.Sin(Time.time * 5f) * 3f : 0, 8f * dt);
            Quaternion trucos = Quaternion.Euler(-mortalAcum + bamboleo, giroAcum + giroVisualVert, inclinacion);
            pivote.localRotation = trucos;
            bici.manubrio.localRotation = Quaternion.Euler(0, direccionVisual + barspin, 0);
            if (ciclista != null)
            {
                Vector3 pos = Vector3.zero; Quaternion rot = Quaternion.identity;
                if (poseActiva)
                {
                    if (poseNombre == "Superman") { pos = new Vector3(0, .25f, -.45f); rot = Quaternion.Euler(-70, 0, 0); }
                    else if (poseNombre == "Sin manos") { pos = new Vector3(0, .18f, -.05f); rot = Quaternion.Euler(-12, 0, 0); }
                    else { pos = new Vector3(.35f, .1f, 0); rot = Quaternion.Euler(0, 0, -28); } // can-can
                }
                ciclista.raiz.localPosition = Vector3.Lerp(ciclista.raiz.localPosition, pos, 14f * dt);
                ciclista.raiz.localRotation = Quaternion.Slerp(ciclista.raiz.localRotation, rot, 14f * dt);
            }
        }
    }
}
