using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cromacorre
{
    /// <summary>
    /// Dónde está la cámara:
    ///  • Tercera persona: detrás y arriba del slime, girando con la gravedad.
    ///  • Primera persona: desde los ojos del slime.
    ///  • Realidad virtual: pantalla dividida (visor tipo cartón) y giroscopio; inclinar la cabeza gira.
    ///  • Realidad aumentada: la cámara del teléfono de fondo y la torre como maqueta delante de ti.
    /// </summary>
    public class Vistas : MonoBehaviour
    {
        public const int CapaFondo = 30;

        Camera cam, ojoI, ojoD, camFondo;
        Transform cabeza;
        GameObject fondoRA;
        RawImage imagenRA;
        WebCamTexture webcam;
        Quaternion calibracion = Quaternion.identity;
        bool hayGiro;
        public Vista Modo { get; private set; } = Vista.Tercera;

        // gestos de cabeza en RV
        bool brazoLateral = true, brazoAbajo = true;

        public void Iniciar(Camera principal)
        {
            cam = principal;
            cabeza = new GameObject("CabezaRV").transform;
            ojoI = CrearOjo("OjoIzquierdo", new Rect(0f, 0f, 0.5f, 1f), -0.032f);
            ojoD = CrearOjo("OjoDerecho", new Rect(0.5f, 0f, 0.5f, 1f), 0.032f);
            cabeza.gameObject.SetActive(false);
        }

        Camera CrearOjo(string nombre, Rect rect, float x)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(cabeza, false);
            go.transform.localPosition = new Vector3(x, 0, 0);
            var c = go.AddComponent<Camera>();
            c.CopyFrom(cam);
            c.rect = rect;
            c.fieldOfView = 80f;
            c.nearClipPlane = 0.03f;
            return c;
        }

        public void Aplicar(Vista v, Transform mundo, Vector3 centroNivel)
        {
            Modo = v;
            bool rv = v == Vista.RV, ra = v == Vista.RA;
            cabeza.gameObject.SetActive(rv);
            cam.enabled = !rv;
            foreach (var ojo in new[] { ojoI, ojoD })
            {
                ojo.clearFlags = CameraClearFlags.Skybox;
                ojo.backgroundColor = cam.backgroundColor;
                ojo.cullingMask = ~(1 << CapaFondo);
            }
            Screen.orientation = rv ? ScreenOrientation.LandscapeLeft : ScreenOrientation.Portrait;

            hayGiro = false;
            if (rv || ra)
            {
                var s = AttitudeSensor.current;
                if (s != null) { InputSystem.EnableDevice(s); hayGiro = true; }
                Calibrar();
            }
            // Realidad aumentada: fondo con la cámara y el mundo como maqueta
            if (ra) EncenderRA(); else ApagarRA();
            if (ra)
            {
                float escala = 0.07f;
                Quaternion yaw = Quaternion.Euler(0, cam.transform.eulerAngles.y, 0);
                cam.transform.position = Vector3.zero;
                mundo.localScale = Vector3.one * escala;
                mundo.rotation = yaw;
                Vector3 ancla = yaw * new Vector3(0, -0.35f, 1.1f);
                mundo.position = ancla - mundo.rotation * (centroNivel * escala);
                cam.clearFlags = CameraClearFlags.Depth;
                cam.cullingMask = ~(1 << CapaFondo);
            }
            else
            {
                mundo.localScale = Vector3.one;
                mundo.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.cullingMask = ~(1 << CapaFondo);
            }
        }

        /// <summary>En RA el mundo sigue al centro del nivel actual.</summary>
        public void RecentrarRA(Transform mundo, Vector3 centroNivel)
        {
            if (Modo != Vista.RA) return;
            Vector3 ancla = mundo.rotation * new Vector3(0, -0.35f, 1.1f);
            mundo.position = ancla - mundo.rotation * (centroNivel * mundo.localScale.x);
        }

        void EncenderRA()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera);
#endif
            if (fondoRA == null)
            {
                var camGO = new GameObject("CamaraFondoRA");
                camFondo = camGO.AddComponent<Camera>();
                camFondo.depth = cam.depth - 1;
                camFondo.clearFlags = CameraClearFlags.SolidColor;
                camFondo.backgroundColor = Color.black;
                camFondo.cullingMask = 1 << CapaFondo;
                fondoRA = new GameObject("FondoRA");
                fondoRA.layer = CapaFondo;
                var canvas = fondoRA.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camFondo;
                canvas.planeDistance = 5f;
                var img = new GameObject("Video");
                img.layer = CapaFondo;
                img.transform.SetParent(fondoRA.transform, false);
                imagenRA = img.AddComponent<RawImage>();
                var r = imagenRA.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            }
            camFondo.gameObject.SetActive(true);
            fondoRA.SetActive(true);
            if (webcam == null && WebCamTexture.devices.Length > 0)
            {
                string nombre = WebCamTexture.devices[0].name;
                foreach (var d in WebCamTexture.devices) if (!d.isFrontFacing) { nombre = d.name; break; }
                webcam = new WebCamTexture(nombre, 1280, 720, 30);
            }
            if (webcam != null) { webcam.Play(); imagenRA.texture = webcam; }
        }

        void ApagarRA()
        {
            if (webcam != null && webcam.isPlaying) webcam.Stop();
            if (fondoRA != null) fondoRA.SetActive(false);
            if (camFondo != null) camFondo.gameObject.SetActive(false);
        }

        Quaternion Giroscopio()
        {
            var s = AttitudeSensor.current;
            if (!hayGiro || s == null) return Quaternion.identity;
            Quaternion q = s.attitude.ReadValue();
            Quaternion r = Quaternion.Euler(90f, 0f, 0f) * new Quaternion(q.x, q.y, -q.z, -q.w);
            if (Screen.orientation == ScreenOrientation.LandscapeLeft) r *= Quaternion.Euler(0, 0, -90f);
            return r;
        }

        public void Calibrar()
        {
            var g = Giroscopio();
            calibracion = Quaternion.Euler(0, -g.eulerAngles.y, 0);
        }

        Quaternion Cabeza => calibracion * Giroscopio();

        /// <summary>Coloca la cámara según el modo. 'corredor' es el slime.</summary>
        public void Seguir(Transform corredor, bool instantaneo)
        {
            if (corredor == null) return;
            Vector3 arriba = corredor.up, frente = corredor.forward;
            float kp = instantaneo ? 1f : 1f - Mathf.Exp(-7f * Time.deltaTime);
            float kr = instantaneo ? 1f : 1f - Mathf.Exp(-6f * Time.deltaTime);
            switch (Modo)
            {
                case Vista.Tercera:
                {
                    Vector3 objetivo = corredor.position + arriba * 1.75f - frente * 3.1f;
                    Quaternion mirar = Quaternion.LookRotation(corredor.position + frente * 1.8f + arriba * 0.2f - objetivo, arriba);
                    cam.transform.position = Vector3.Lerp(cam.transform.position, objetivo, kp);
                    cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, mirar, kr);
                    cam.fieldOfView = 62f;
                    break;
                }
                case Vista.Primera:
                {
                    Vector3 objetivo = corredor.position + arriba * 0.12f + frente * 0.05f;
                    Quaternion mirar = Quaternion.LookRotation(frente * 3f - arriba * 0.6f, arriba);
                    cam.transform.position = objetivo;
                    cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, mirar, instantaneo ? 1f : 1f - Mathf.Exp(-12f * Time.deltaTime));
                    cam.fieldOfView = 78f;
                    break;
                }
                case Vista.RV:
                {
                    cabeza.position = corredor.position + arriba * 0.15f;
                    Quaternion baseRot = Quaternion.LookRotation(frente, arriba);
                    cabeza.rotation = Quaternion.Slerp(cabeza.rotation, baseRot * Cabeza, instantaneo ? 1f : 1f - Mathf.Exp(-15f * Time.deltaTime));
                    cam.transform.SetPositionAndRotation(cabeza.position, cabeza.rotation);
                    break;
                }
                case Vista.RA:
                {
                    cam.transform.position = Vector3.zero;
                    cam.transform.rotation = hayGiro ? Cabeza : Quaternion.Euler(30f, 0, 0);
                    cam.fieldOfView = 60f;
                    AjustarVideo();
                    break;
                }
            }
        }

        void AjustarVideo()
        {
            if (webcam == null || imagenRA == null || webcam.width < 32) return;
            var r = imagenRA.rectTransform;
            var canvas = (RectTransform)fondoRA.transform;
            float giro = -webcam.videoRotationAngle;
            bool rotada = Mathf.Abs(webcam.videoRotationAngle) % 180 != 0;
            float w = webcam.width, h = webcam.height;
            float cw = canvas.rect.width, ch = canvas.rect.height;
            float ancho = rotada ? h : w, alto = rotada ? w : h;
            float escala = Mathf.Max(cw / ancho, ch / alto);
            r.sizeDelta = new Vector2(w * escala, h * escala);
            r.localEulerAngles = new Vector3(0, 0, giro);
            r.localScale = new Vector3(1f, webcam.videoVerticallyMirrored ? -1f : 1f, 1f);
        }

        /// <summary>Gestos de cabeza en RV: inclinar a un lado gira; mirar abajo pasa por debajo.</summary>
        public Entrada GestoCabeza()
        {
            if (Modo != Vista.RV || !hayGiro) return Entrada.Ninguna;
            Vector3 e = Cabeza.eulerAngles;
            float roll = Mathf.DeltaAngle(0, e.z), pitch = Mathf.DeltaAngle(0, e.x);
            Entrada r = Entrada.Ninguna;
            if (Mathf.Abs(roll) < 10f) brazoLateral = true;
            else if (brazoLateral && Mathf.Abs(roll) > 22f) { brazoLateral = false; r = roll > 0 ? Entrada.Izquierda : Entrada.Derecha; }
            if (pitch < 12f) brazoAbajo = true;
            else if (brazoAbajo && pitch > 30f) { brazoAbajo = false; r = Entrada.Abajo; }
            return r;
        }

        public void Apagar()
        {
            ApagarRA();
            Screen.orientation = ScreenOrientation.Portrait;
        }

        public static string Nombre(Vista v)
        {
            switch (v)
            {
                case Vista.Primera: return "1ª persona";
                case Vista.RV: return "Realidad virtual";
                case Vista.RA: return "Realidad aumentada";
                default: return "3ª persona";
            }
        }
    }
}
