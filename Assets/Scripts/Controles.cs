using UnityEngine;

namespace PedalExpress
{
    /// <summary>
    /// Controles táctiles (multitoque) y de teclado.
    /// Izquierda: palanca virtual (girar; abajo = frenar; arriba = pedalear si el autopedaleo está apagado).
    /// Derecha: SALTO (mantén para cargar), y según el momento GIRO / MORTAL / POSE (en el aire) o MANUAL (en el suelo).
    /// Teclado: WASD o flechas, Espacio salto, J giro, K mortal, L pose, Shift manual, B timbre, Esc pausa, M mapa.
    /// </summary>
    public static class Controles
    {
        public static float Giro, Pedal;
        public static bool Salto, Truco360, Mortal, Pose, Manual, Habilitado = true, AutoPedal = true;
        public static bool SaltoSoltado, Timbre, Pausa, Mapa, Telefono;
        public static Vector2 PalancaCentro, PalancaPos;
        public static bool PalancaActiva;

        static int dedoPalanca = -1;

        // Botones (en coordenadas GUI: origen arriba a la izquierda, píxeles)
        public static Rect BotonSalto, BotonGiro, BotonMortal, BotonPose, BotonManual, BotonTimbre;

        public static void Distribuir()
        {
            float u = Mathf.Min(Screen.width, Screen.height) / 6.2f;
            float W = Screen.width, H = Screen.height;
            BotonSalto = new Rect(W - u * 1.55f, H - u * 1.55f, u * 1.35f, u * 1.35f);
            BotonGiro = new Rect(W - u * 2.75f, H - u * 1.25f, u, u);
            BotonMortal = new Rect(W - u * 2.45f, H - u * 2.45f, u, u);
            BotonPose = new Rect(W - u * 1.3f, H - u * 2.75f, u, u);
            BotonManual = BotonGiro;
            BotonTimbre = new Rect(W - u * .8f, H * .42f, u * .65f, u * .65f);
        }

        static bool En(Rect r, Vector2 gui) => (gui - r.center).magnitude < r.width * .58f;

        public static void Actualizar()
        {
            Distribuir();
            bool saltoAntes = Salto;
            Giro = 0; Pedal = AutoPedal ? 1f : 0f;
            Salto = Truco360 = Mortal = Pose = Manual = false;
            Timbre = Pausa = Mapa = Telefono = false;
            PalancaActiva = false;
            if (!Habilitado) { dedoPalanca = -1; SaltoSoltado = false; return; }

            // ---------------------------------------------------------- táctil
            bool dedoVivo = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                Vector2 gui = new Vector2(t.position.x, Screen.height - t.position.y);
                bool termina = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                if (t.phase == TouchPhase.Began && dedoPalanca < 0 && gui.x < Screen.width * .45f && gui.y > Screen.height * .3f)
                {
                    dedoPalanca = t.fingerId;
                    PalancaCentro = gui;
                }
                if (t.fingerId == dedoPalanca)
                {
                    if (termina) { dedoPalanca = -1; continue; }
                    dedoVivo = true;
                    float radio = Mathf.Min(Screen.width, Screen.height) * .12f;
                    Vector2 d = (gui - PalancaCentro) / radio;
                    if (d.magnitude > 1) { PalancaCentro += (gui - PalancaCentro) - (gui - PalancaCentro).normalized * radio; d = d.normalized; }
                    PalancaPos = gui;
                    PalancaActiva = true;
                    Giro = Mathf.Abs(d.x) < .12f ? 0 : d.x;
                    float y = -d.y; // arriba positivo
                    if (y < -.35f) Pedal = Mathf.Lerp(0, -1, (-y - .35f) / .65f);
                    else if (!AutoPedal) Pedal = Mathf.Clamp01(y * 1.5f);
                    continue;
                }
                if (termina) continue;
                if (En(BotonSalto, gui)) Salto = true;
                else if (En(BotonGiro, gui)) { Truco360 = true; Manual = true; }
                else if (En(BotonMortal, gui)) Mortal = true;
                else if (En(BotonPose, gui)) Pose = true;
                else if (t.phase == TouchPhase.Began && En(BotonTimbre, gui)) Timbre = true;
            }
            if (!dedoVivo) dedoPalanca = -1;

            // ---------------------------------------------------------- teclado
            float h = 0, v = 0;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1;
            if (h != 0) Giro = h;
            if (v < 0) Pedal = -1;
            else if (v > 0) Pedal = 1;
            if (Input.GetKey(KeyCode.Space)) Salto = true;
            if (Input.GetKey(KeyCode.J)) Truco360 = true;
            if (Input.GetKey(KeyCode.K)) Mortal = true;
            if (Input.GetKey(KeyCode.L)) Pose = true;
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) Manual = true;
            if (Input.GetKeyDown(KeyCode.B)) Timbre = true;
            if (Input.GetKeyDown(KeyCode.Escape)) Pausa = true;
            if (Input.GetKeyDown(KeyCode.M)) Mapa = true;
            if (Input.GetKeyDown(KeyCode.P)) Telefono = true;

            if (saltoAntes && !Salto) SaltoSoltado = true; // se consume en FixedUpdate
        }
    }
}
