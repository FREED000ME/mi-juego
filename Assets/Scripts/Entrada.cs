using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chatarra
{
    public enum Maniobra { Ninguna, TonelI, TonelD, Rizo, Picada }
    public enum ModoVuelo { Planeo, Directo, Joystick }

    /// <summary>Tamaño de pantalla y unidad dp. Las pruebas lo fijan a mano.</summary>
    public static class Pantalla
    {
        public static int fijoW, fijoH; public static float fijoU;
        public static float W { get { return fijoW > 0 ? fijoW : Screen.width; } }
        public static float H { get { return fijoH > 0 ? fijoH : Screen.height; } }
        public static float U
        {
            get
            {
                if (fijoU > 0) return fijoU;
                float u = Screen.dpi > 60 ? Screen.dpi / 160f : H / 380f;
                return Mathf.Clamp(u, H / 480f, H / 330f);
            }
        }
        public static Rect Segura { get { return fijoW > 0 ? new Rect(0, 0, fijoW, fijoH) : Screen.safeArea; } }
    }

    /// <summary>
    /// Inclinación del teléfono + gestos de los pulgares.
    /// La inclinación se mide contra la gravedad (sensor que Android calcula con giroscopio y acelerómetro):
    /// no deriva y funciona sentado o acostado.
    /// </summary>
    public class Entrada
    {
        public Vector2 eje; public float gas = .6f;
        public bool fuego, especial, escudo, turbo, pulso, cambiarArma, pausa; public Maniobra maniobra;
        public float frote; public bool haySensor; public string sensor = "";
        public System.Action<Entrada, float> piloto; // piloto automático para las pruebas

        Vector3 grav = Vector3.down, neutra = Vector3.down; float sinSenal, discrepa;
        Vector2 ejeSuave;

        class Dedo { public int id; public Vector2 ini, pos, ant; public float t; public string rol; public bool usado; public float gasIni; public readonly List<Vector3> h = new List<Vector3>(); }
        readonly List<Dedo> dedos = new List<Dedo>();
        float ultimoToqueIzq = -9, pellizcoHasta;

        // ---------------------------------------------------------------- posiciones de los controles, en dp
        static float Izq { get { return Pantalla.Segura.xMin / Pantalla.U; } }
        static float Der { get { return Pantalla.Segura.xMax / Pantalla.U; } }
        static float Aba { get { return Pantalla.Segura.yMin / Pantalla.U; } }
        static float Arr { get { return Pantalla.Segura.yMax / Pantalla.U; } }
        public static Vector3 BFuego { get { return new Vector3(Der - 88, Aba + 84, 46); } }
        public static Vector3 BEspecial { get { return new Vector3(Der - 186, Aba + 62, 34); } }
        public static Vector3 BArma { get { return new Vector3(Der - 66, Aba + 188, 32); } }
        public static Vector3 BEscudo { get { return new Vector3(Izq + 156, Aba + 62, 34); } }
        public static Vector3 BPausa { get { return new Vector3(Der - 44, Arr - 40, 20); } }
        public static Vector3 BCentrar { get { return new Vector3(Izq + 44, Arr - 40, 20); } }
        public static Rect Gas { get { return new Rect(Izq + 42, Aba + 48, 34, 170); } }
        static bool En(Vector2 p, Vector3 b, float extra = 1.2f) { return (p - (Vector2)b).magnitude < b.z * extra; }

        // ---------------------------------------------------------------- sensor
        public void ActivarSensor()
        {
            if (GravitySensor.current != null) { InputSystem.EnableDevice(GravitySensor.current); sensor = "giroscopio"; haySensor = true; }
            else if (SystemInfo.supportsAccelerometer) { sensor = "acelerómetro"; haySensor = true; }
            else { sensor = "joystick"; haySensor = false; }
            Input.compensateSensors = true;
        }
        void LeerSensor(float dt)
        {
            Vector3 g = Vector3.zero, ac = Input.acceleration;
            if (GravitySensor.current != null && sinSenal < .6f) g = GravitySensor.current.gravity.ReadValue();
            if (g.sqrMagnitude < .01f)
            {
                sinSenal += dt; g = Input.acceleration;
                if (g.sqrMagnitude < .01f) return;
                grav = Vector3.Slerp(grav, g.normalized, 1 - Mathf.Exp(-dt * 9)); return;
            }
            // si el sensor de gravedad contradice al acelerómetro en reposo, se confía en el acelerómetro
            if (Mathf.Abs(ac.magnitude - 1) < .15f) { discrepa = Mathf.Max(0, discrepa + (Vector3.Dot(g.normalized, ac.normalized) < .6f ? dt : -dt)); if (discrepa > 1) sinSenal = 99; }
            grav = Vector3.Slerp(grav, g.normalized, 1 - Mathf.Exp(-dt / .06f));
        }
        public void Centrar() { neutra = grav; ejeSuave = Vector2.zero; }
        static float Alabeo(Vector3 g) { return Mathf.Asin(Mathf.Clamp(g.x, -1, 1)) * Mathf.Rad2Deg; }
        static float Cabeceo(Vector3 g) { return Mathf.Atan2(-g.y, -g.z) * Mathf.Rad2Deg; }
        static float Curva(float grados, float max)
        {
            float a = Mathf.Clamp01((Mathf.Abs(grados) - 2) / (max - 2));
            return Mathf.Sign(grados) * Mathf.Pow(a, 1.4f);
        }

        /// <summary>Paso intermedio de un cuadro lento: lo sostenido sigue, los toques no se repiten.</summary>
        public void SoloMantener() { turbo = pulso = cambiarArma = pausa = false; maniobra = Maniobra.Ninguna; frote = 0; }
        // ---------------------------------------------------------------- cada cuadro
        public void Tick(float dt)
        {
            turbo = pulso = cambiarArma = pausa = false; maniobra = Maniobra.Ninguna; frote = 0;
            if (piloto != null) { piloto(this, dt); return; }
            LeerSensor(dt);
            var op = Juego.I.op;
            Vector2 e = Vector2.zero;
            if (op.modo != ModoVuelo.Joystick && haySensor)
            {
                float max = Mathf.Lerp(34, 16, op.sensibilidad);
                e.x = Curva(Alabeo(grav) - Alabeo(neutra), max);
                e.y = Curva(Mathf.DeltaAngle(Cabeceo(neutra), Cabeceo(grav)), max * .85f) * (op.invertir ? -1 : 1);
            }
            Tocar(ref e, op);
            Teclado(ref e);
            ejeSuave = Vector2.Lerp(ejeSuave, e, 1 - Mathf.Exp(-dt / .05f));
            eje = Vector2.ClampMagnitude(ejeSuave, 1.15f);
        }

        void Tocar(ref Vector2 e, Opciones op)
        {
            float u = Pantalla.U, ahora = Time.unscaledTime, medio = Pantalla.W / u * .42f;
            fuego = op.autofuego; especial = false; bool escudoBoton = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i); Vector2 p = t.position / u;
                var d = dedos.Find(x => x.id == t.fingerId);
                if (t.phase == UnityEngine.TouchPhase.Began)
                {
                    if (d != null) dedos.Remove(d);
                    d = new Dedo { id = t.fingerId, ini = p, pos = p, ant = p, t = ahora, gasIni = gas, rol = Rol(p, medio) };
                    dedos.Add(d);
                    if (d.rol == "pausa") pausa = true;
                    if (d.rol == "centrar") { Centrar(); Juego.I.ui.Aviso("CENTRADO"); Vibrar.Corto(); }
                    if (d.rol == "arma") cambiarArma = true;
                    if (d.rol == "gas") { if (ahora - ultimoToqueIzq < .32f) { turbo = true; ultimoToqueIzq = -9; } else ultimoToqueIzq = ahora; }
                }
                if (d == null) continue;
                d.ant = d.pos; d.pos = p; d.h.Add(new Vector3(p.x, p.y, ahora));
                while (d.h.Count > 2 && ahora - d.h[0].z > .30f) d.h.RemoveAt(0);
                if (t.phase == UnityEngine.TouchPhase.Ended || t.phase == UnityEngine.TouchPhase.Canceled) { Deslizar(d, ahora); dedos.Remove(d); }
            }
            if (Input.touchCount == 0) dedos.Clear();

            Dedo iz = null, de = null;
            foreach (var d in dedos)
            {
                if (d.ini.x < medio) iz = d; else de = d;
                if (d.rol == "fuego") fuego = true;
                if (d.rol == "especial") especial = true;
                if (d.rol == "escudo") escudoBoton = true;
                if (d.rol == "gas")
                {
                    if (op.modo == ModoVuelo.Joystick || !haySensor) { e = Vector2.ClampMagnitude((d.pos - d.ini) / 55f, 1); gas = .68f; }
                    else gas = Mathf.Clamp01(d.gasIni + (d.pos.y - d.ini.y) / 130f);
                }
                if (d.rol == "libre" || d.rol == "gas") frote += Mathf.Abs(d.pos.x - d.ant.x);
            }
            // dos pulgares: juntar = escudo, separar = pulso. La defensa siempre gana.
            if (iz != null && de != null)
            {
                float a = iz.pos.x - iz.h[0].x, b = de.pos.x - de.h[0].x;
                if (a > 32 && b < -32) { pellizcoHasta = float.MaxValue; iz.usado = de.usado = true; }
                else if (a < -32 && b > 32 && !iz.usado && !de.usado) { pulso = true; iz.usado = de.usado = true; }
            }
            else pellizcoHasta = 0;
            escudo = escudoBoton || pellizcoHasta > ahora;
            foreach (var d in dedos) Deslizar(d, ahora);
        }
        static string Rol(Vector2 p, float medio)
        {
            if (En(p, BPausa, 1.5f)) return "pausa";
            if (En(p, BCentrar, 1.5f)) return "centrar";
            if (En(p, BFuego)) return "fuego";
            if (En(p, BEspecial)) return "especial";
            if (En(p, BArma)) return "arma";
            if (En(p, BEscudo)) return "escudo";
            return p.x < medio ? "gas" : "libre";
        }
        /// <summary>60 dp en menos de 200 ms con el pulgar derecho.</summary>
        void Deslizar(Dedo d, float ahora)
        {
            if (d.usado || (d.rol != "libre" && d.rol != "fuego")) return;
            Vector2 desde = d.pos; foreach (var q in d.h) if (ahora - q.z <= .2f) { desde = q; break; }
            Vector2 v = d.pos - desde; if (v.magnitude < 60) return;
            // si el otro pulgar viene al encuentro, puede ser un pellizco: se espera
            foreach (var o in dedos) if (o != d && o.h.Count > 1 && (o.pos.x - o.h[0].x) * v.x < -12 * Mathf.Abs(v.x) && Mathf.Abs(v.x) > Mathf.Abs(v.y)) return;
            d.usado = true;
            if (Mathf.Abs(v.x) > Mathf.Abs(v.y)) maniobra = v.x < 0 ? Maniobra.TonelI : Maniobra.TonelD;
            else maniobra = v.y > 0 ? Maniobra.Rizo : Maniobra.Picada;
        }

        void Teclado(ref Vector2 e)
        {
            if (Application.isMobilePlatform) return;
            e.x += (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
            e.y += (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
            fuego |= Input.GetKey(KeyCode.Space); especial |= Input.GetKey(KeyCode.F); escudo |= Input.GetKey(KeyCode.LeftShift);
            if (Input.GetKeyDown(KeyCode.Tab)) cambiarArma = true;
            if (Input.GetKeyDown(KeyCode.Q)) maniobra = Maniobra.TonelI;
            if (Input.GetKeyDown(KeyCode.E)) maniobra = Maniobra.TonelD;
            if (Input.GetKeyDown(KeyCode.R)) maniobra = Maniobra.Rizo;
            if (Input.GetKeyDown(KeyCode.C)) maniobra = Maniobra.Picada;
            if (Input.GetKeyDown(KeyCode.X)) pulso = true;
            if (Input.GetKeyDown(KeyCode.T)) turbo = true;
            gas = Mathf.Clamp01(gas + Input.mouseScrollDelta.y * .1f);
        }
        public void Reiniciar() { dedos.Clear(); gas = .6f; pellizcoHasta = 0; fuego = especial = escudo = false; eje = ejeSuave = Vector2.zero; }
    }

    public static class Vibrar
    {
        public static void Corto() { Ms(18, 90); }
        public static void Golpe() { Ms(70, 220); }
        public static void Ms(long ms, int fuerza)
        {
            if (Juego.I == null || !Juego.I.op.vibrar || Application.platform != RuntimePlatform.Android) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (vib == null)
                {
                    using (var v = new AndroidJavaClass("android.os.Build$VERSION")) api = v.GetStatic<int>("SDK_INT");
                    using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var act = up.GetStatic<AndroidJavaObject>("currentActivity")) vib = act.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                if (api >= 26)
                {
                    using (var ef = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var e = ef.CallStatic<AndroidJavaObject>("createOneShot", ms, fuerza)) vib.Call("vibrate", e);
                }
                else vib.Call("vibrate", ms);
            }
            catch (System.Exception) { if (ms > 60) Handheld.Vibrate(); }
#endif
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vib; static int api;
#endif
    }
}
