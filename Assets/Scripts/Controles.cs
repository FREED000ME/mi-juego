using System.Collections.Generic;
using UnityEngine;

namespace PedalExpress
{
    public enum Gesto { Arriba, Abajo, Izquierda, Derecha, Pellizcar, Abrir, DosDedos }

    /// <summary>
    /// Controles de Pedal Express.
    /// • Dos botones: PEDAL IZQUIERDO y PEDAL DERECHO. Hay que alternarlos para avanzar: más ritmo = más velocidad.
    ///   Mantener los dos a la vez = frenar.
    /// • Giroscopio: inclina el teléfono como volante para girar; un movimiento brusco hacia arriba = salto.
    /// • Pantalla táctil (fuera de los pedales), en el aire: deslizar arriba = mortal atrás, abajo = mortal adelante,
    ///   izquierda/derecha = giro 360, pellizcar = sin manos, abrir dos dedos = Superman, toque con dos dedos = barspin,
    ///   mantener un dedo = can-can. En el suelo: deslizar arriba/abajo = manual.
    /// • Modo "botones" (ajustes o teléfonos sin sensores): palanca para girar y botón de salto.
    /// • Teclado (editor): Z/X pedales (alternar), A/D girar, Espacio saltar, flechas = gestos, Q pellizcar, E abrir,
    ///   R dos dedos, F mantener, B timbre, Esc pausa, M mapa, P pedidos, Tab mochila.
    /// </summary>
    public static class Controles
    {
        public static float Giro, Pedal, Cadencia;
        public static bool Freno, Habilitado = true, Manteniendo;
        public static bool Timbre, Pausa, Mapa, Telefono, Mochila;
        public static bool ModoBotones;          // palanca + botón de salto en lugar de sensores
        public static bool InvertirGiro;
        public static float Sensibilidad = 1f;   // 0.5 .. 2
        public static float SaltoFuerza;         // >0 cuando hay un salto pendiente (0..1)
        public static readonly Queue<Gesto> Gestos = new Queue<Gesto>();
        public static int UltimoPedal;           // -1 izq, 1 der (para animar las piernas)
        public static float InclinacionVista;    // grados, para dibujar el volante
        public static bool HaySensor => SystemInfo.supportsAccelerometer;

        // Botones en píxeles (origen arriba a la izquierda)
        public static Rect PedalIzq, PedalDer, BotonSalto, BotonTimbre, BotonCentrar;
        public static Vector2 PalancaCentro, PalancaPos;
        public static bool PalancaActiva, PedalIzqPresionado, PedalDerPresionado;

        static readonly List<float> golpes = new List<float>();
        static int ladoAnterior;
        static float calibracion, enfriarSalto, filtroY;
        static Vector3 accBaja;
        static int dedoPalanca = -1;
        static bool sensoresListos;
        static float ambosDesde = -1f;

        class Dedo { public Vector2 inicio; public float t0; public bool usado, enBoton; }
        static readonly Dictionary<int, Dedo> dedos = new Dictionary<int, Dedo>();
        static float distPellizco = -1f;
        static bool pellizcoUsado;

        public static void Distribuir()
        {
            float W = Screen.width, H = Screen.height, u = Mathf.Min(W, H) / 5.2f;
            PedalIzq = new Rect(u * .25f, H - u * 1.45f, u * 1.2f, u * 1.2f);
            PedalDer = new Rect(W - u * 1.45f, H - u * 1.45f, u * 1.2f, u * 1.2f);
            BotonSalto = new Rect(W - u * 2.75f, H - u * 1.2f, u * .95f, u * .95f);
            BotonTimbre = new Rect(W - u * .8f, H * .42f, u * .6f, u * .6f);
            BotonCentrar = new Rect(u * .25f, H * .42f, u * .6f, u * .6f);
        }

        static bool En(Rect r, Vector2 gui) => (gui - r.center).magnitude < r.width * .62f;

        public static void Centrar() { calibracion = AnguloSensor(); }

        static float AnguloSensor()
        {
            // Con Input.compensateSensors (activado) la aceleración ya viene en ejes de la pantalla:
            // x = derecha de la pantalla, y = arriba de la pantalla, z = hacia afuera.
            // El volante es el giro del teléfono dentro del plano de la pantalla (como un volante de auto);
            // inclinarlo hacia adelante o atrás no cambia este ángulo.
            Vector3 a = Input.acceleration;
            Vector2 g = new Vector2(a.x, a.y);
            if (g.magnitude < .2f) return calibracion;
            return Mathf.Atan2(g.x, -g.y) * Mathf.Rad2Deg;
        }

        public static void Actualizar()
        {
            Distribuir();
            if (!sensoresListos)
            {
                sensoresListos = true;
                Input.compensateSensors = true;
                if (SystemInfo.supportsGyroscope) Input.gyro.enabled = true;
                accBaja = Input.acceleration;
            }
            float ahora = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            Giro = 0; Freno = false; Manteniendo = false;
            Timbre = Pausa = Mapa = Telefono = Mochila = false;
            PalancaActiva = PedalIzqPresionado = PedalDerPresionado = false;
            if (!Habilitado) { dedos.Clear(); dedoPalanca = -1; Gestos.Clear(); SaltoFuerza = 0; golpes.Clear(); Pedal = Cadencia = 0; return; }

            // ------------------------------------------------------------ táctil
            int tocandoPantalla = 0;
            var libres = new List<Touch>();
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                Vector2 gui = new Vector2(t.position.x, Screen.height - t.position.y);
                bool termina = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                if (t.phase == TouchPhase.Began)
                {
                    var d = new Dedo { inicio = gui, t0 = ahora };
                    if (En(PedalIzq, gui)) { Golpe(-1, ahora); d.enBoton = true; }
                    else if (En(PedalDer, gui)) { Golpe(1, ahora); d.enBoton = true; }
                    else if (En(BotonTimbre, gui)) { Timbre = true; d.enBoton = true; }
                    else if (En(BotonCentrar, gui)) { Centrar(); d.enBoton = true; }
                    else if (ModoBotones && En(BotonSalto, gui)) { SaltoFuerza = .7f; d.enBoton = true; }
                    else if (ModoBotones && dedoPalanca < 0 && gui.x < Screen.width * .45f && gui.y > Screen.height * .25f && gui.y < Screen.height - Mathf.Min(Screen.width, Screen.height) / 5.2f * 1.6f)
                    { dedoPalanca = t.fingerId; PalancaCentro = gui; d.enBoton = true; }
                    dedos[t.fingerId] = d;
                }
                if (!dedos.TryGetValue(t.fingerId, out var dedo)) { dedo = new Dedo { inicio = gui, t0 = ahora }; dedos[t.fingerId] = dedo; }

                if (En(PedalIzq, gui) && !termina) PedalIzqPresionado = true;
                if (En(PedalDer, gui) && !termina) PedalDerPresionado = true;

                if (t.fingerId == dedoPalanca)
                {
                    if (termina) { dedoPalanca = -1; }
                    else
                    {
                        float radio = Mathf.Min(Screen.width, Screen.height) * .11f;
                        Vector2 dd = (gui - PalancaCentro) / radio;
                        if (dd.magnitude > 1) { PalancaCentro = gui - (gui - PalancaCentro).normalized * radio; dd = dd.normalized; }
                        PalancaPos = gui; PalancaActiva = true;
                        Giro = Mathf.Abs(dd.x) < .1f ? 0 : dd.x;
                    }
                }
                else if (!dedo.enBoton)
                {
                    if (!termina) { tocandoPantalla++; libres.Add(t); }
                    Vector2 mov = gui - dedo.inicio;
                    float umbral = Mathf.Max(40f, Screen.dpi > 0 ? Screen.dpi * .25f : 60f);
                    if (!dedo.usado && mov.magnitude > umbral && Input.touchCount == 1)
                    {
                        dedo.usado = true;
                        if (Mathf.Abs(mov.y) > Mathf.Abs(mov.x)) Gestos.Enqueue(mov.y < 0 ? Gesto.Arriba : Gesto.Abajo);
                        else Gestos.Enqueue(mov.x > 0 ? Gesto.Derecha : Gesto.Izquierda);
                    }
                    if (!termina && !dedo.usado && Input.touchCount == 1 && ahora - dedo.t0 > .4f && mov.magnitude < umbral * .6f) Manteniendo = true;
                }
                if (termina) dedos.Remove(t.fingerId);
            }

            // dos dedos: pellizcar, abrir o tocar
            if (libres.Count == 2)
            {
                float dist = Vector2.Distance(libres[0].position, libres[1].position);
                if (distPellizco < 0) { distPellizco = dist; pellizcoUsado = false; }
                else if (!pellizcoUsado)
                {
                    if (dist < distPellizco * .65f) { Gestos.Enqueue(Gesto.Pellizcar); pellizcoUsado = true; Marcar(libres); }
                    else if (dist > distPellizco * 1.5f) { Gestos.Enqueue(Gesto.Abrir); pellizcoUsado = true; Marcar(libres); }
                }
            }
            else if (distPellizco >= 0)
            {
                // toque rápido con dos dedos que no se movieron
                if (!pellizcoUsado && libres.Count < 2) Gestos.Enqueue(Gesto.DosDedos);
                distPellizco = -1f;
            }

            // ------------------------------------------------------------ sensores
            if (!ModoBotones && HaySensor && dedoPalanca < 0)
            {
                float ang = Mathf.DeltaAngle(calibracion, AnguloSensor());
                InclinacionVista = Mathf.Lerp(InclinacionVista, ang, 12f * dt);
                float g = InclinacionVista / 30f * Sensibilidad;
                if (Mathf.Abs(InclinacionVista) < 3.5f) g = 0;
                Giro = Mathf.Clamp(InvertirGiro ? -g : g, -1f, 1f);

                // salto: aceleración brusca hacia arriba o giro rápido del teléfono hacia arriba
                enfriarSalto -= dt;
                float subida = 0;
                if (SystemInfo.supportsGyroscope && Input.gyro.enabled)
                {
                    Vector3 grav = Input.gyro.gravity;
                    if (grav.sqrMagnitude > .01f) subida = -Vector3.Dot(Input.gyro.userAcceleration, grav.normalized);
                    // tirón del teléfono hacia ti (giro rápido sobre el eje horizontal de la pantalla)
                    float cabeceo = Mathf.Abs(Input.gyro.rotationRateUnbiased.x);
                    if (cabeceo > 6f) subida = Mathf.Max(subida, .6f + (cabeceo - 6f) * .12f);
                }
                else
                {
                    Vector3 a = Input.acceleration;
                    accBaja = Vector3.Lerp(accBaja, a, 3f * dt);
                    Vector3 alta = a - accBaja;
                    subida = -Vector3.Dot(alta, accBaja.normalized);
                }
                filtroY = Mathf.Max(subida, filtroY - dt * 3f);
                if (enfriarSalto <= 0 && subida > .55f)
                {
                    SaltoFuerza = Mathf.Clamp01((subida - .55f) / .9f) * .7f + .3f;
                    enfriarSalto = .6f;
                }
            }

            // ------------------------------------------------------------ teclado (editor y pruebas)
            if (Input.GetKeyDown(KeyCode.Z)) Golpe(-1, ahora);
            if (Input.GetKeyDown(KeyCode.X)) Golpe(1, ahora);
            if (Input.GetKey(KeyCode.Z) && Input.GetKey(KeyCode.X)) { PedalIzqPresionado = PedalDerPresionado = true; }
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) && !Input.GetKey(KeyCode.LeftShift)) Giro = -1;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) && !Input.GetKey(KeyCode.LeftShift)) Giro = 1;
            if (Input.GetKeyDown(KeyCode.Space)) SaltoFuerza = .8f;
            if (Input.GetKey(KeyCode.LeftShift))
            {
                if (Input.GetKeyDown(KeyCode.UpArrow)) Gestos.Enqueue(Gesto.Arriba);
                if (Input.GetKeyDown(KeyCode.DownArrow)) Gestos.Enqueue(Gesto.Abajo);
                if (Input.GetKeyDown(KeyCode.LeftArrow)) Gestos.Enqueue(Gesto.Izquierda);
                if (Input.GetKeyDown(KeyCode.RightArrow)) Gestos.Enqueue(Gesto.Derecha);
            }
            if (Input.GetKeyDown(KeyCode.Q)) Gestos.Enqueue(Gesto.Pellizcar);
            if (Input.GetKeyDown(KeyCode.E)) Gestos.Enqueue(Gesto.Abrir);
            if (Input.GetKeyDown(KeyCode.R)) Gestos.Enqueue(Gesto.DosDedos);
            if (Input.GetKey(KeyCode.F)) Manteniendo = true;
            if (Input.GetKeyDown(KeyCode.B)) Timbre = true;
            if (Input.GetKeyDown(KeyCode.Escape)) Pausa = true;
            if (Input.GetKeyDown(KeyCode.M)) Mapa = true;
            if (Input.GetKeyDown(KeyCode.P)) Telefono = true;
            if (Input.GetKeyDown(KeyCode.Tab)) Mochila = true;
            if (Input.GetKeyDown(KeyCode.C)) Centrar();
            if (Gestos.Count > 6) Gestos.Dequeue();

            // ------------------------------------------------------------ ritmo de pedaleo
            if (PedalIzqPresionado && PedalDerPresionado)
            {
                if (ambosDesde < 0) ambosDesde = ahora;
                if (ahora - ambosDesde > .15f) Freno = true;
            }
            else ambosDesde = -1f;
            golpes.RemoveAll(x => ahora - x > 1.4f);
            float suma = 0;
            foreach (var g in golpes) suma += 1f;
            Cadencia = Mathf.Lerp(Cadencia, suma / 1.4f, 6f * dt);            // golpes por segundo efectivos
            float objetivo = Freno ? 0 : Mathf.Clamp01(Cadencia / 3.6f);     // ~3.6 pedaladas por segundo = fuerza total
            Pedal = Mathf.MoveTowards(Pedal, objetivo, dt * (objetivo > Pedal ? 6f : 1.6f));
        }

        static void Marcar(List<Touch> ts)
        {
            foreach (var t in ts) if (dedos.TryGetValue(t.fingerId, out var d)) d.usado = true;
        }

        /// <summary>Un pedalazo. Alternar izquierda y derecha cuenta completo; repetir el mismo lado cuenta 30 %.</summary>
        static void Golpe(int lado, float ahora)
        {
            bool alterna = lado != ladoAnterior;
            if (alterna) golpes.Add(ahora);
            else if (golpes.Count == 0 || ahora - golpes[golpes.Count - 1] > .2f) { golpes.Add(ahora); if (golpes.Count > 1 && Random.value > .3f) golpes.RemoveAt(golpes.Count - 1); }
            ladoAnterior = lado;
            UltimoPedal = lado;
        }

        public static bool SacarGesto(out Gesto g)
        {
            if (Gestos.Count > 0) { g = Gestos.Dequeue(); return true; }
            g = Gesto.Arriba; return false;
        }
    }
}
